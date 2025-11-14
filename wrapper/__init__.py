"""
BioGaze Wrapper Package
Wrapper Python para integração do BioGaze com outras aplicações
"""

from .biogaze_wrapper import avaliar_imagem, inicializar, obter_features, BioGazeEvaluator

__all__ = ['avaliar_imagem', 'inicializar', 'obter_features', 'BioGazeEvaluator']
